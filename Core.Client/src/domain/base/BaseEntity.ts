import IBaseEntity from '../interfaces/IBaseEntity'

export abstract class BaseEntity implements IBaseEntity {
    id: string

    constructor(id: string) {
        this.id = id
    }
}

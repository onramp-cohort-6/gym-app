import IBaseEntity from './IBaseEntity'

export default interface IAuditableEntity extends IBaseEntity {
    createdAt: string
    createdBy: string
    lastModifiedAt: string | null
    lastModifiedBy: string | null
}
